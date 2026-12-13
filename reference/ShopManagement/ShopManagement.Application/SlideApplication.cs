using _0_Framework.Application;
using ShopManagement.Application.Contracts.Slide;
using ShopManagement.Domain.SlideAgg;

namespace ShopManagement.Application
{
    public class SlideApplication : ISlideApplication
    {
        #region constractor
         readonly ISlideRepository _slideRepository;
         readonly IFileUploader _fileUploader;

        public SlideApplication(ISlideRepository slideRepository, IFileUploader fileUploader)
        {
            _slideRepository = slideRepository;
            _fileUploader = fileUploader;
        }
        #endregion

        #region create slide
        public OperationResult CreateSlide(CreateSlide command)
        {
            var operation = new OperationResult();
            var pictureName = _fileUploader.Upload(command.Picture, "Slides");
            var slide = new Slide(pictureName, command.PictureAlt, command.PictureTitle,
                command.Heading, command.Title, command.Text, command.BtnText, command.Link);
            _slideRepository.Create(slide);
            _slideRepository.SaveChanges();
            return operation.Succedded();
        }
        #endregion

        #region edit slide
        public OperationResult EditSlide(EditSlide command)
        {
            var operation = new OperationResult();
            var slide = _slideRepository.GetById(command.Id);
            if (slide == null)
                return operation.Failed(ApplicationMessages.RecordNotFound, NotificationType.Warning);

            var pictureName = _fileUploader.Upload(command.Picture, "Slides");
            slide.Edit(pictureName, command.PictureAlt, command.PictureTitle, command.Heading,
                command.Title, command.Text, command.BtnText, command.Link);
            _slideRepository.SaveChanges();
            return operation.Succedded("عملیات ویرایش اسلاید با موفقیت انجام شد");

        }
        #endregion

        #region get slide details
        public EditSlide GetDetails(long id)
        {
            return _slideRepository.GetDetails(id);
        }
        #endregion

        #region get slide list
        public List<SlideViewModel> GetSlideList()
        {
            return _slideRepository.GetSlideList();
        }
        #endregion

        #region remove slide
        public OperationResult RemoveSlide(long id)
        {
            var operation = new OperationResult();
            var slide = _slideRepository.GetById(id);
            if (slide == null)
                return operation.Failed(ApplicationMessages.RecordNotFound);

            slide.Remove();
            _slideRepository.SaveChanges();
            return operation.Succedded("عملیات حذف اسلاید با موفقیت انجام شد");
        }
        #endregion

        #region restore slide
        public OperationResult RestoreSlide(long id)
        {
            var operation = new OperationResult();
            var slide = _slideRepository.GetById(id);
            if (slide == null)
                return operation.Failed(ApplicationMessages.RecordNotFound);

            slide.Restore();
            _slideRepository.SaveChanges();
            return operation.Succedded("عملیات بازگردانی اسلاید با موفقیت انجام شد");
        }
        #endregion

    }
}
